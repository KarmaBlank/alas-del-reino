// Traducido de test/features/mount/bird_status_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;


/// <summary>Con una roca de 3 u.</summary>
public partial class RockWorld : FakeWorld
{
    public Vector3 Rock;

    public override Vector3 ObstaclePush(Vector3 p, double radius)
    {
        var c = Rock;
        if ((c is null) || p.DistanceTo(c) > radius + 3L)
        {
            return null;
        }
        return p.Normalized();
    }
}

/// <summary>Del tamaño del planeta: mar de un lado y lomas del otro.</summary>
public partial class BigWorld : FakeWorld
{
    public const double R = 12500.0;

    public override bool IsWater(Vector3 d)
    {
        return d.X < 0L;
    }

    public override double SurfaceRadius(Vector3 d)
    {
        return IsWater(d) ? R + 500L : R + 20L * (D.Mod((d.X * 300L), 1L));
    }
}
public static partial class BirdStatusTestLib
{
    public const double _dt = 0.008333333333333333;
    public static readonly BirdGenome _genome = BirdGenome.FromSeed(3L);

    public static RideState _near(double? birdZ = default)
    {
        var rider = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + 0.12, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        // Al lado: su cuerpo a 0,4 u (`mount.md` §15.7).
        var birdPos = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, birdZ ?? (0.8 * BirdStatusTestLib._genome.BodyRadius + 0.4)).Normalized();
        var bird = new BirdState(genome: BirdStatusTestLib._genome, body: new FlightState(position: birdPos * (FlightPhysicsTestLib.RadiusOf + 1L + BirdStatusTestLib._genome.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0)));
        return new RideState(rider: rider, bird: bird);
    }

    public static void _run(Ride ride, RideState r, double seconds, FlightInput input = null)
    {
        input ??= FlightInput.None;
        for (long i = 0; i < seconds * 120L; i++)
        {
            ride.Step(r, input, BirdStatusTestLib._dt);
        }
    }

    /// <summary>`mount.md` §16: el ave salvaje, domada o descansando.</summary>
    public static void MainOf()
    {
        Comprobar.Test("por defecto es tuya (partidas viejas y --medir)", () => { Comprobar.Expect(BirdStatusTestLib._near().Status, BirdStatus.Tame); });
        Comprobar.Test("salvaje: no se monta, no viene con la X ni con la E", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            r.Status = BirdStatus.Wild;
            r.Nest = r.Bird.Body.Position.Clone();
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsFalse);
            ride.Call(r);
            Comprobar.Expect(r.Bird.Mode, Comprobar.IsNot(BirdMode.Coming));
            BirdStatusTestLib._run(ride, r, 0.5, new FlightInput(interact: true));
            Comprobar.Expect(r.Mounted || r.Mounting, Comprobar.IsFalse);
            Comprobar.Expect(r.Status, BirdStatus.Wild);
        });
        Comprobar.Test("salvaje: cerca se puede domar; ya domada se monta", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            r.Status = BirdStatus.Wild;
            BirdStatusTestLib._run(ride, r, 0.2);
            Comprobar.Expect(ride.CanTame(r), Comprobar.IsTrue);
            ride.Tame(r);
            Comprobar.Expect(r.Status, BirdStatus.Tame);
            Comprobar.Expect(ride.CanTame(r), Comprobar.IsFalse);
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsTrue);
        });
        Comprobar.Test("salvaje lejos: no se puede domar", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near(birdZ: 20.0);
            r.Status = BirdStatus.Wild;
            Comprobar.Expect(ride.CanTame(r), Comprobar.IsFalse);
        });
        Comprobar.Test("salvaje apartada vuelve a su nido", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near(birdZ: 8.0);
            r.Status = BirdStatus.Wild;
            var nestDir = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 2.0).Normalized();
            r.Nest = nestDir * (FlightPhysicsTestLib.RadiusOf + 1L + BirdStatusTestLib._genome.GroundOffset);
            BirdStatusTestLib._run(ride, r, 8.0);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(r.Nest), Comprobar.LessThan(1L));
        });
        Comprobar.Test("descansando: se va, desaparece y no te atrapa", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            ride.Rest(r);
            Comprobar.Expect(r.Status, BirdStatus.Resting);
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsFalse);
            BirdStatusTestLib._run(ride, r, Ride.RestFade + 0.1);
            Comprobar.Expect(Ride.Hidden(r), Comprobar.IsTrue);
            Comprobar.Expect(Ride.Fade(r), 0L);
            // E no la llama ni la monta.
            BirdStatusTestLib._run(ride, r, 0.2, new FlightInput(interact: true));
            Comprobar.Expect(r.Status, BirdStatus.Resting);
        });
        Comprobar.Test("descansando: la X la vuelve tuya y viene", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            ride.Rest(r);
            BirdStatusTestLib._run(ride, r, Ride.RestFade + 0.1);
            ride.Call(r);
            Comprobar.Expect(r.Status, BirdStatus.Tame);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Coming);
            Comprobar.Expect(Ride.Hidden(r), Comprobar.IsFalse);
        });
        Comprobar.Test("montada no se va a descansar", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            ride.MountNow(r);
            ride.Rest(r);
            Comprobar.Expect(r.Status, BirdStatus.Tame);
        });
        Comprobar.Test("el nido: igual con la misma semilla y sobre el suelo", () =>
        {
            var world = new FakeWorld();
            var start = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L, 0.0);
            var a = Ride.NestFor(world, start, 42L, 0.5);
            var b = Ride.NestFor(world, start, 42L, 0.5);
            var c = Ride.NestFor(world, start, 43L, 0.5);
            Comprobar.Expect(a, b);
            Comprobar.Expect(a, Comprobar.IsNot(c));
            Comprobar.Expect(a.Length, Comprobar.CloseTo(FlightPhysicsTestLib.RadiusOf + 1L + 0.5, 1e-3));
        });
        Comprobar.Test("el nido queda a 300–700 u, en la cima y nunca en el agua", () =>
        {
            var world = new BigWorld();
            var start = Vector3.Create(0.0, BigWorld.R, 0.0);
            for (long s = 0; s < 10; s++)
            {
                double d = Ride.NestFor(world, start, s, 0.5).DistanceTo(start);
                Comprobar.Expect(d, Comprobar.InInclusiveRange(Ride.NestMin * 0.9, Ride.NestMax * 1.02));
                Comprobar.Expect(world.IsWater(Ride.NestFor(world, start, s, 0.5).Normalized()), Comprobar.IsFalse);
            }
        });
        Comprobar.Test("si la cima tiene una roca, el nido se corre al claro", () =>
        {
            var world = new RockWorld();
            var ride = new Ride(world: world, genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near(birdZ: 20.0);
            r.Status = BirdStatus.Wild;
            r.Nest = r.Bird.Body.Position.Clone();
            world.Rock = r.Nest.Clone();
            BirdStatusTestLib._run(ride, r, 15.0);
            Comprobar.Expect(r.Nest.DistanceTo(world.Rock), Comprobar.GreaterThan(Ride.NestClear));
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(r.Nest), Comprobar.LessThan(1.5));
        });
        Comprobar.Test("en la prueba se monta pero no es tuya hasta el final", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            r.Status = BirdStatus.Wild;
            r.Nest = r.Bird.Body.Position.Clone();
            Comprobar.Expect(ride.TryWild(r), Comprobar.IsTrue);
            BirdStatusTestLib._run(ride, r, 1.0);
            Comprobar.Expect(r.Mounted, Comprobar.IsTrue);
            Comprobar.Expect(r.Status, BirdStatus.Wild);
            ride.EndWild(r, tamed: true);
            Comprobar.Expect(r.Mounted, Comprobar.IsTrue);
            Comprobar.Expect(r.Status, BirdStatus.Tame);
        });
        Comprobar.Test("si te tira, ruedas y vuelve a su nido", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near();
            r.Status = BirdStatus.Wild;
            r.Nest = r.Bird.Body.Position.Clone();
            ride.TryWild(r);
            BirdStatusTestLib._run(ride, r, 1.0);
            ride.EndWild(r, tamed: false, thrown: true);
            Comprobar.Expect(r.Mounted, Comprobar.IsFalse);
            Comprobar.Expect(r.Rider.Tumble, Comprobar.GreaterThan(0L));
            Comprobar.Expect(r.Status, BirdStatus.Wild);
            BirdStatusTestLib._run(ride, r, 10.0);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(r.Nest), Comprobar.LessThan(1.5));
        });
        Comprobar.Test("de lejos se la ve dar vueltas sobre su cima", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStatusTestLib._genome);
            var r = BirdStatusTestLib._near(birdZ: 100.0);
            r.Status = BirdStatus.Wild;
            r.Nest = r.Bird.Body.Position.Clone();
            double ground = r.Nest.Length;
            BirdStatusTestLib._run(ride, r, Ride.NestCycle - 5L);
            Comprobar.Expect(r.Bird.Body.Position.Length - ground, Comprobar.GreaterThan(15L));
            BirdStatusTestLib._run(ride, r, 25.0);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(r.Nest), Comprobar.LessThan(1.5));
        });
        Comprobar.Test("copiar conserva el estado y el nido", () =>
        {
            var r = BirdStatusTestLib._near();
            r.Status = BirdStatus.Wild;
            r.Nest = Vector3.Create(1.0, 2.0, 3.0);
            var c = r.Copy();
            Comprobar.Expect(c.Status, BirdStatus.Wild);
            Comprobar.Expect(c.Nest, Vector3.Create(1.0, 2.0, 3.0));
        });
    }
}
