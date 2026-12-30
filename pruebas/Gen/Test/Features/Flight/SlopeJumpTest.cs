// Traducido de test/features/flight/slope_jump_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>Una ladera recta que sube [k] u por cada u hacia +z.</summary>
public partial class SlopeJumpTestSlope : FakeWorld
{
    public readonly double K;

    public SlopeJumpTestSlope(double k)
    {
        this.K = k;
    }

    public override double SurfaceRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + 1L + K * d.Z * FlightPhysicsTestLib.RadiusOf;
    }

    public override double FloorRadius(Vector3 d)
    {
        return SurfaceRadius(d);
    }
}
public static partial class SlopeJumpTestLib
{

    /// <summary>
    /// Lo más que se aleja del suelo de debajo al saltar (u), quieta o
    /// corriendo hacia +z.
    /// </summary>
    public static double _jump(FlightTuning t, double k, bool run)
    {
        var p = new FlightPhysics(world: new SlopeJumpTestSlope(k), canFly: false, tuning: t);
        var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + t.GroundOffset, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0));
        const double dt = 0.008333333333333333;
        FlightInput input(bool jump = false)
        {
            return new FlightInput(walk: run ? (Vector3)(s.Forward.Clone()) : (Vector3)(null), action: jump);
        }
        for (long i = 0; i < 360; i++)
        {
            p.Step(s, input(), dt);
        }
        double peak = 0.0;
        for (long i = 0; i < 240; i++)
        {
            p.Step(s, input(jump: i < 20), dt);
            var d = s.Position.Normalized();
            double air = s.Position.Length - p.World.SurfaceRadius(d) - t.GroundOffset;
            if (air > peak)
            {
                peak = air;
            }
        }
        return peak;
    }

    /// <summary>
    /// Saltar corriendo cuesta arriba (`criaturas.md` §4.3.2): lo que subía
    /// por la cuesta se conserva al despegar.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test(("montada: corriendo, en el llano y cuesta arriba, salta como " + "quieta"), () =>
        {
            foreach (long n in DartList<long>.Of(new long[] { 40L, 46L, 21L }))
            {
                var t = MountTuning.ForGenome(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(n), 1L));
                double still = SlopeJumpTestLib._jump(t, 0.0, run: false);
                Comprobar.Expect(still, Comprobar.GreaterThan(1L), reason: $"#{n}");
                foreach (double k in DartList<double>.Of(new double[] { 0.0, 0.4, 0.7 }))
                {
                    double run = SlopeJumpTestLib._jump(t, k, run: true);
                    Comprobar.Expect(run, Comprobar.GreaterThan(0.95 * still), reason: $"#{n} cuesta {D.S(k)}");
                    // Sin salir disparada: como mucho un 35 % más.
                    Comprobar.Expect(run, Comprobar.LessThan(1.35 * still), reason: $"#{n} cuesta {D.S(k)}");
                }
            }
        });
        Comprobar.Test("a pie, cuesta abajo el salto no se acorta por la cuesta", () =>
        {
            var t = FlightTuning.Traveler;
            double flat = SlopeJumpTestLib._jump(t, 0.0, run: true);
            Comprobar.Expect(SlopeJumpTestLib._jump(t, -0.4, run: true), Comprobar.GreaterThan(0.9 * flat));
        });
    }
}
