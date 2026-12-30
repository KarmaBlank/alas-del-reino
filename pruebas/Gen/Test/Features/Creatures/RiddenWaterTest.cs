// Traducido de test/features/creatures/ridden_water_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Una montura de agua montada en mar hondo (10 u): la física del jinete
/// y el cuerpo llevado como en `CreatureController._carry` (resorte a la
/// silla con lo vertical, salto bajo el jinete a más de 3 u y la cara
/// hacia donde mira el jinete).
/// </summary>
public partial class Ridden
{
    public readonly CreatureGenome G;
    public readonly FlightTuning Tuning;
    public FlightPhysics Physics;
    public FlightState Rider;
    public CreatureBody Body;

    public Ridden(SpeciesDef s)
    {
        this.G = CreatureGenome.Create(s, 1L);
        this.Tuning = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
        Physics = new FlightPhysics(world: new FakeWorld(ground: -10.0), tuning: Tuning, canFly: false);
        var o1_ = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + Tuning.GroundOffset, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0));
        o1_.InWater = true;
        Rider = o1_;
        double seat = MountTuning.SaddleHeight(G);
        Body = new CreatureBody(G, position: Rider.Position - Vector3.Create(0.0, seat, 0.0), ground: new LocalGround(point: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf - 10L, 0.0), waterHeight: 10.0));
        // Que se acomode bajo el jinete.
        for (long i = 0; i < 120; i++)
        {
            Carry();
            Body.Step(RiddenWaterTestLib._dt);
        }
    }

    public double Seat
    {
        get => MountTuning.SaddleHeight(G);
    }

    /// <summary>Lo que falta para que la silla quede bajo el jinete (u).</summary>
    public Vector3 Gap
    {
        get
        {
            var up = Rider.Position.Normalized();
            return (Rider.Position - (up * Seat)) - Body.SaddleSpine;
        }
    }

    public void Carry()
    {
        var up = Rider.Position.Normalized();
        var err = Gap;
        if (err.Length > 3L)
        {
            Body.Teleport(Body.Center + err);
            return;
        }
        var fwd = Rider.Forward - (up * Rider.Forward.Dot(up));
        if (fwd.Length2 > 1e-8)
        {
            fwd.Normalize();
        }
        var o2_ = Body;
        o2_.Ridden = true;
        o2_.DesiredVelocity.SetFrom(Rider.Velocity + (err * 6.0));
        o2_.FaceTarget = Body.Center + (Rider.Forward * 10.0);
        o2_.LookTarget = Body.HeadPosition + (fwd * 5.0);
    }

    public void Step(FlightInput input)
    {
        Physics.Step(Rider, input, RiddenWaterTestLib._dt);
        Carry();
        Body.Step(RiddenWaterTestLib._dt);
    }
}
public static partial class RiddenWaterTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// `criaturas.md` §7.3.8: montada en el agua no gira sola y, con C,
    /// bucea con el jinete.
    /// </summary>
    public static void MainOf()
    {
        var water = D.Build(new DartList<SpeciesDef>(), l3_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.Rideable && (s.Mount == MountKind.Water))
                {
                    l3_.Add(s);
                }
            }
        });
        Comprobar.Test("hay acuáticas montables y las anfibias no bucean", () =>
        {
            Comprobar.Expect(water, Comprobar.IsNotEmpty);
            foreach (var s in CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s2) => s2.Mount == MountKind.Amphibious))
            {
                Comprobar.Expect(MountTuning.ForGenome(CreatureGenome.Create(s, 1L)).SurfaceDive, Comprobar.IsFalse, reason: s.Name);
            }
        });
        foreach (var s in water)
        {
            Comprobar.Test($"{s.Name}: montada y sin tocar nada, 30 s quieta", () =>
            {
                var r = new Ridden(s);
                var f0 = r.Body.Forward.Clone();
                var r0 = r.Rider.Forward.Clone();
                double worst = 0.0;
                for (long i = 0; i < 30L * 60L; i++)
                {
                    r.Step(new FlightInput());
                    var f = r.Body.Forward;
                    worst = System.Math.Max(worst, System.Math.Acos(D.Clamp((double)f.Dot(f0), -1.0, 1.0)));
                }
                double riderTurn = System.Math.Acos(D.Clamp((double)r.Rider.Forward.Dot(r0), -1.0, 1.0));
                Comprobar.Expect(riderTurn, Comprobar.LessThan((5L * System.Math.PI) / 180L), reason: s.Name);
                Comprobar.Expect(worst, Comprobar.LessThan((5L * System.Math.PI) / 180L), reason: s.Name);
            });
            Comprobar.Test($"{s.Name}: montado, C bucea con la criatura", () =>
            {
                var r = new Ridden(s);
                double top0 = r.Rider.Position.Length;
                double worstGap = 0.0;
                for (long i = 0; i < 4L * 60L; i++)
                {
                    r.Step(new FlightInput(descend: true));
                    worstGap = System.Math.Max(worstGap, r.Gap.Length);
                }
                Comprobar.Expect(r.Rider.Mode, MotionMode.Diving, reason: s.Name);
                Comprobar.Expect(top0 - r.Rider.Position.Length, Comprobar.GreaterThan(0.8), reason: s.Name);
                // La criatura baja con él todo el tiempo: lo dibujado del jinete va
                // a su silla y se corre a lo más 0,6 × tamaño (`_seatRider`).
                Comprobar.Expect(worstGap, Comprobar.LessThan(0.6 * r.G.Size), reason: s.Name);
            });
        }
    }
}
