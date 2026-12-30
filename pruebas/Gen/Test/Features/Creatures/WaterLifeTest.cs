// Traducido de test/features/creatures/water_life_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>Tierra en x &lt; 2 u del polo; mar de 5 u de hondo del otro lado.</summary>
public partial class WaterLifeTestShore : FakeWorld
{

    public WaterLifeTestShore()
    {
    }

    public static bool _sea(Vector3 d)
    {
        return d.X * FlightPhysicsTestLib.RadiusOf > 2L;
    }

    public override double SurfaceRadius(Vector3 d)
    {
        return _sea(d) ? FlightPhysicsTestLib.RadiusOf : FlightPhysicsTestLib.RadiusOf + 1L;
    }

    public override double FloorRadius(Vector3 d)
    {
        return _sea(d) ? FlightPhysicsTestLib.RadiusOf - 5L : FlightPhysicsTestLib.RadiusOf + 1L;
    }

    public override bool IsWater(Vector3 d)
    {
        return _sea(d);
    }
}
public static partial class WaterLifeTestLib
{
    public static readonly BirdGenome _bird = BirdGenome.FromSeed(3L);

    /// <summary>`mount.md` §18 y `criaturas.md` §18.</summary>
    public static void MainOf()
    {
        Comprobar.Group("El ave no se para en el agua (mount.md §18)", () =>
        {
            Comprobar.Test("busca tierra cerca; sin tierra, nada", () =>
            {
                var pilot = new BirdPilot(new WaterLifeTestShore());
                var overSea = Vector3.Create(5.0, FlightPhysicsTestLib.RadiusOf, 0.0).Normalized() * FlightPhysicsTestLib.RadiusOf;
                var dry = pilot.DryNear(overSea, 0.2);
                Comprobar.Expect(WaterLifeTestShore._sea(dry.Normalized()), Comprobar.IsFalse);
                Comprobar.Expect(dry.DistanceTo(overSea), Comprobar.LessThan(15L));
                var open = new BirdPilot(new FakeWorld(ground: -5.0));
                Comprobar.Expect(open.DryNear(Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 0.0), 0.2), Comprobar.IsNull);
            });
            Comprobar.Test("sola sobre el agua queda suspendida, sin bajar a ella", () =>
            {
                var ride = new Ride(world: new WaterLifeTestShore(), genome: WaterLifeTestLib._bird);
                var dir = Vector3.Create(6.0, FlightPhysicsTestLib.RadiusOf, 0.0).Normalized();
                var r = new RideState(rider: new FlightState(position: Vector3.Create(-1.0, FlightPhysicsTestLib.RadiusOf + 1.12, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0)), bird: new BirdState(genome: WaterLifeTestLib._bird, body: new FlightState(position: dir * (FlightPhysicsTestLib.RadiusOf + 1L), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Airborne)));
                ride.Pilot.Settle(r.Bird);
                Comprobar.Expect(r.Bird.Body.IsGrounded, Comprobar.IsFalse);
                double lowest = DartDouble.Infinity;
                for (long i = 0; i < 120L * 5L; i++)
                {
                    ride.Step(r, FlightInput.None, (double)1L / 120L);
                    var b = r.Bird.Body;
                    Comprobar.Expect(b.IsGrounded, Comprobar.IsFalse);
                    lowest = System.Math.Min(lowest, b.Position.Length - FlightPhysicsTestLib.RadiusOf - WaterLifeTestLib._bird.GroundOffset);
                }
                Comprobar.Expect(lowest, Comprobar.GreaterThan(BirdPilot.HoverLift(WaterLifeTestLib._bird.Size) - 0.3));
            });
            Comprobar.Test("montada, baja despacio al agua y la roza sin posarse", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: -5.0), tuning: WaterLifeTestLib._bird.Tuning);
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1.5, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Airborne, speed: 4.0);
                for (long i = 0; i < 60L * 6L; i++)
                {
                    p.Step(s, FlightInput.None, (double)1L / 60L);
                    Comprobar.Expect(s.IsGrounded, Comprobar.IsFalse);
                    Comprobar.Expect(s.Position.Length, Comprobar.GreaterThanOrEqualTo(FlightPhysicsTestLib.RadiusOf + WaterLifeTestLib._bird.GroundOffset - 1e-6));
                }
            });
        });
        Comprobar.Group("Montura de agua: bucear con C (mount.md §18.4)", () =>
        {
            var water = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Mount == MountKind.Water));
            var land = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Mount == MountKind.Land));
            FlightState swim(double offset)
            {
                var o1_ = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + offset, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0));
                o1_.InWater = true;
                return o1_;
            }
            Comprobar.Test("C en la superficie bucea solo en las de agua", () =>
            {
                var t = MountTuning.ForGenome(CreatureGenome.Create(water, 2L));
                Comprobar.Expect(t.SurfaceDive, Comprobar.IsTrue);
                var p = new FlightPhysics(world: new FakeWorld(ground: -10.0), tuning: t, canFly: false);
                var s = swim(t.GroundOffset);
                for (long i = 0; i < 30; i++)
                {
                    p.Step(s, new FlightInput(descend: true), (double)1L / 60L);
                }
                Comprobar.Expect(s.Mode, MotionMode.Diving);
                Comprobar.Expect(s.Position.Length, Comprobar.LessThan(FlightPhysicsTestLib.RadiusOf));
                var tl = MountTuning.ForGenome(CreatureGenome.Create(land, 2L));
                var pl = new FlightPhysics(world: new FakeWorld(ground: -10.0), tuning: tl, canFly: false);
                var sl = swim(tl.GroundOffset);
                for (long i = 0; i < 30; i++)
                {
                    pl.Step(sl, new FlightInput(descend: true), (double)1L / 60L);
                }
                Comprobar.Expect(sl.Mode, MotionMode.Grounded);
            });
        });
        Comprobar.Group("Criaturas y agua (criaturas.md §18)", () =>
        {
            var walker = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Plan == BodyPlan.Quadruped) && (!s.Aquatic) && (s.LegCount == 4));
            double midHeight(CreatureBody b)
            {
                var m = b.Spine.Point(D.DivInt(b.Spine.Count, 2));
                return b.Ground.HeightOf(m.X, m.Y, m.Z);
            }
            Comprobar.Test("en agua honda flota con el lomo a ras y no se hunde", () =>
            {
                var g = CreatureGenome.Create(walker, 5L);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround(waterHeight: 6.0));
                for (long i = 0; i < 60L * 10L; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, (i < 300) ? 1.0 : 0.0);
                    b.Step((double)1L / 60L);
                }
                Comprobar.Expect(b.Swimming, Comprobar.IsTrue);
                double r = b.Spine.Radii[D.DivInt(b.Spine.Count, 2)];
                Comprobar.Expect(midHeight(b), Comprobar.CloseTo(6L - r * CreatureBody.FloatSink, System.Math.Max(r * 0.6, 0.1)));
            });
            Comprobar.Test("en agua baja camina por el fondo", () =>
            {
                var g = CreatureGenome.Create(walker, 5L);
                var dry = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                var wet = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround(waterHeight: 0.05));
                for (long i = 0; i < 60L * 3L; i++)
                {
                    dry.Step((double)1L / 60L);
                    wet.Step((double)1L / 60L);
                }
                Comprobar.Expect(wet.Swimming, Comprobar.IsFalse);
                Comprobar.Expect(midHeight(wet), Comprobar.CloseTo(midHeight(dry), 0.02));
            });
            Comprobar.Test("al pasear evita el agua", () =>
            {
                double maxX(System.Func<Vector3, bool> avoid = null)
                {
                    var brain = new CreatureBrain(temperament: Temperament.Curious, active: ActiveTime.Always, home: new Vector3(default(Vector3.CtorZero)), size: 1.0, seed: 11L);
                    brain.Avoid = avoid;
                    var p = new Vector3(default(Vector3.CtorZero));
                    double most = 0.0;
                    for (long i = 0; i < 10L * 400L; i++)
                    {
                        brain.Decide(0.1, p, Vector3.Create(0.0, 0.0, 1.0), new DartList<PlayerSighting>());
                        p.AddScaled(brain.DesiredVelocity, 0.1);
                        most = System.Math.Max(most, p.X);
                    }
                    return most;
                }
                Comprobar.Expect(maxX(), Comprobar.GreaterThan(5L));
                // sin evitar, cruza
                Comprobar.Expect(maxX(avoid: (Vector3 p) => p.X > 2L), Comprobar.LessThan(2.5));
            });
            Comprobar.Test("la nadadora en nado de superficie sube hasta el jinete", () =>
            {
                // La nadadora más grande (en una chica la diferencia no se ve).
                var fish = ((SpeciesDef)(object)(D.Also(CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && s.Aquatic && ((s.Plan == BodyPlan.Fish) || (s.Plan == BodyPlan.Manta) || (s.Plan == BodyPlan.Serpent))).ToList(), o2_ => { o2_.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(b.MaxSize, a.MaxSize)); })).First);
                double top(bool surface)
                {
                    var b = new CreatureBody(CreatureGenome.Create(fish, 3L), position: Vector3.Create(0.0, 8.0, 0.0), ground: new LocalGround(waterHeight: 10.0));
                    b.SurfaceSwim = surface;
                    for (long i = 0; i < 60L * 15L; i++)
                    {
                        var h = b.HeadPosition;
                        b.DesiredVelocity.SetValues(1.0, D.Clamp((double)(9.95 - h.Y), -1.0, 1.0), 0.0);
                        b.Step((double)1L / 60L);
                    }
                    return b.HeadPosition.Y;
                }
                double r = new CreatureBody(CreatureGenome.Create(fish, 3L), position: new Vector3(default(Vector3.CtorZero))).Spine.Radii[0];
                Comprobar.Expect(top(surface: false), Comprobar.LessThanOrEqualTo(10L - r * 1.5 + 0.05));
                Comprobar.Expect(top(surface: true), Comprobar.GreaterThan(10L - r * 1.5 + 0.1));
            });
        });
    }
}
