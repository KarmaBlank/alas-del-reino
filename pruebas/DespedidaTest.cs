#nullable disable
using Worldloom.Features.Coop.Domain;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Mount.Domain;
using Worldloom.Test.Features.Mount;
namespace Worldloom.Test.Features.Creatures;

/// <summary>Despedir y llamar con su cuerpo (`criaturas.md` §7.1.1).</summary>
public static class DespedidaTestLib
{
    const double R = 1000.0, Dt = 1.0 / 60.0;
    static readonly Vector3 Me = Vector3.Create(0.0, R, 0.0);
    static Vector3 On(double x, double z) => Vector3.Create(x, R, z).Normalized() * R;

    /// <summary>Camina la despedida [s] segundos a [speed]; devuelve dónde quedó.</summary>
    static Vector3 Walk(Parting p, Vector3 at, double s, double speed, System.Func<Vector3, bool> open, System.Action<Vector3> each = null)
    {
        for (long i = 0; i < s / Dt; i++)
        {
            p.Step(Dt, at, open);
            if (p.Heading is not null) at = (at + p.Heading * (speed * Dt)).Normalized() * R;
            each?.Invoke(at);
        }
        return at;
    }

    public static void MainOf()
    {
        Comprobar.Test("se aleja de ti y se funde con la distancia, sin volver a verse", () =>
        {
            var p = new Parting(PartingWay.Walk, Me, On(2, 0), 1.0);
            double last = 1.0;
            p.Step(Dt, On(2, 0), _ => true);
            Comprobar.Expect(p.Shown, 1.0);
            var end = Walk(p, On(2, 0), 6.0, 3.0, _ => true, at =>
            {
                if (at.DistanceTo(On(2, 0)) < 6.5) Comprobar.Expect(p.Shown, 1.0);
                Comprobar.Expect(p.Shown <= last, true);
                last = p.Shown;
            });
            Comprobar.Expect(p.Shown, 0.0);
            Comprobar.Expect(end.X > 16.0 && System.Math.Abs(end.Z) < 0.5, true, reason: $"{end.X} {end.Z}");
        });
        Comprobar.Test("encerrada, se queda quieta y se funde igual", () =>
        {
            var p = new Parting(PartingWay.Walk, Me, On(2, 0), 1.0);
            Walk(p, On(2, 0), 6.0, 3.0, _ => false);
            Comprobar.Expect(p.Heading is null, true);
            Comprobar.Expect(p.Shown, 1.0);
            Walk(p, On(2, 0), 3.1, 3.0, _ => false);
            Comprobar.Expect(p.Shown, 0.0);
        });
        Comprobar.Test("la de tierra rodea el agua; la que vuela no pregunta", () =>
        {
            // Un lago delante de ella.
            bool dry(Vector3 q) => q.X < 6.0;
            var p = new Parting(PartingWay.Walk, Me, On(2, 0), 1.0);
            var end = Walk(p, On(2, 0), 8.0, 3.0, dry, at => Comprobar.Expect(dry(at), true));
            Comprobar.Expect(end.DistanceTo(On(2, 0)) > 8.0, true);
            var f = new Parting(PartingWay.Fly, Me, On(2, 0), 1.0);
            Comprobar.Expect(Walk(f, On(2, 0), 3.0, 5.0, dry).X > 12.0, true);
        });
        Comprobar.Test("cómo se va cada una", () =>
        {
            foreach (var s in CreatureFamilyLib.ClassicSpecies)
            {
                var way = Parting.WayOf(s, false);
                Comprobar.Expect(way, CreatureFlight.CanFly(s) ? PartingWay.Fly : s.Aquatic ? PartingWay.Swim : PartingWay.Walk, reason: s.Name);
                double speed = Parting.Speed(way, 1.0, 1.5, 6.0);
                // Alcanza a perderse de vista antes de que se acabe el tiempo.
                Comprobar.Expect(speed * Parting.FadeAfter > 16.0, true, reason: s.Name);
            }
            Comprobar.Expect(Parting.WayOf(CreatureFamilyLib.ClassicSpecies.FirstWhere((SpeciesDef s) => !s.Aquatic && !s.Wings), true), PartingWay.Swim);
        });
        Comprobar.Test("la que llamas entra detrás de lo que ves y con camino", () =>
        {
            var look = Vector3.Create(0.0, 0.0, 1.0);
            var to = On(0, 2);
            var from = SummonPath.From(to, Me, look, SummonPath.Far, _ => true);
            Comprobar.Expect(from.Z < 0.0, true);
            Comprobar.Expect(System.Math.Abs(from.DistanceTo(Me) - 14.0) < 0.2, true);
            // Con una pared a la derecha entra por el otro lado, y nunca la cruza.
            bool open(Vector3 q) => q.X * from.X <= 1.0;
            var other = SummonPath.From(to, Me, look, SummonPath.Far, open);
            Comprobar.Expect(other.X * from.X < 0.0, true);
            Comprobar.Expect(SummonPath.From(to, Me, look, SummonPath.Far, _ => false) is null, true);
            Comprobar.Expect(SummonPath.From(to, Me, look, SummonPath.Close, _ => true).DistanceTo(Me) < 7.2, true);
        });
        Comprobar.Test("el ave: se va volando, se funde lejos y vuelve por detrás", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStoreTestLib._genome);
            var r = BirdStoreTestLib._scene();
            ride.Rest(r);
            BirdStoreTestLib._run(ride, r, 3.0);
            Comprobar.Expect(Ride.Fade(r), 1.0);
            BirdStoreTestLib._run(ride, r, 3.1);
            Comprobar.Expect(Ride.Hidden(r), true);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(r.Rider.Position) > 80.0, true, reason: $"{r.Bird.Body.Position.DistanceTo(r.Rider.Position)}");
            var look = Vector3.Create(1.0, 0.0, 0.0);
            ride.Call(r, look);
            Comprobar.Expect((r.Bird.Body.Position - r.Rider.Position).Dot(look) < -20.0, true);
            Comprobar.Expect(Ride.Fade(r), 0.0);
            BirdStoreTestLib._run(ride, r, 2.0);
            Comprobar.Expect(Ride.Fade(r), 1.0);
            BirdStoreTestLib._run(ride, r, 12.0);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(r.Rider.Position) < 6.0, true, reason: $"{r.Bird.Body.Position.DistanceTo(r.Rider.Position)}");
        });
        Comprobar.Test("cayendo, el ave que descansaba llega a atraparte", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStoreTestLib._genome);
            var r = BirdStoreTestLib._scene();
            ride.Rest(r);
            BirdStoreTestLib._run(ride, r, Ride.RestFade + 0.1);
            r.Rider.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 61L, 0.0);
            r.Rider.Mode = MotionMode.Falling;
            r.Rider.Speed = 6.0;
            ride.Call(r, Vector3.Create(1.0, 0.0, 0.0));
            double t = 0.0;
            while (!r.Mounted && t < 6.0) { ride.Step(r, FlightInput.None, BirdStoreTestLib._dt); t += BirdStoreTestLib._dt; }
            Comprobar.Expect(r.Mounted, true);
            Comprobar.Expect(t < 1.6, true, reason: $"{t}");
        });
        Comprobar.Test("en la sala: la que viene de lejos llega con su lugar, y el ave que descansa se sabe", () =>
        {
            foreach (double far in new[] { 3.0, 14.0, 40.0 })
            {
                var c = CompanionSnapshot.Decode(new CompanionSnapshot(species: 34L, seed: 9L, mode: 2L, dx: far, dy: -1.0, dz: -far, heading: 0.5).Encode());
                Comprobar.Expect(c.Mode, 2L);
                Comprobar.Expect(System.Math.Abs(c.Dx - far) <= 0.26 && System.Math.Abs(c.Dz + far) <= 0.26, true, reason: $"{c.Dx}");
            }
            var r = BirdStoreTestLib._scene();
            var into = BirdStoreTestLib._scene();
            PlayerSnapshot.Decode(PlayerSnapshot.Encode(1L, 1L, 0.0, r), into);
            Comprobar.Expect(into.Status, BirdStatus.Tame);
            r.Status = BirdStatus.Resting;
            r.Bird.Timer = Ride.RestFade;
            PlayerSnapshot.Decode(PlayerSnapshot.Encode(1L, 1L, 0.0, r), into);
            Comprobar.Expect(into.Status, BirdStatus.Resting);
        });
    }
}
