// Traducido de test/features/creatures/mount_weight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MountWeightTestLib
{

    /// <summary>
    /// `criaturas.md` §7.3.4: montada en una terrestre, el andar es firme y
    /// con peso: arranca, frena y gira según el tamaño, traza curvas a toda
    /// carrera y la esquiva es un salto lateral que no la da vuelta.
    /// </summary>
    public static void MainOf()
    {
        const double dt = 0.008333333333333333;
        (FlightPhysics P, FlightState S) rider(CreatureGenome g)
        {
            var t = MountTuning.ForGenome(g);
            var p = new FlightPhysics(world: new FakeWorld(), abilities: BirdLib.WalkerAbilities, tuning: t, canFly: false);
            var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
            return (P: p, S: s);
        }
        // Segundos hasta el 90 % del sprint.
        double timeToSprint(CreatureGenome g)
        {
            (FlightPhysics P, FlightState S) r = rider(g);
            double top = r.P.Tuning.RunSpeed;
            for (long i = 0; i < 1200; i++)
            {
                r.P.Step(r.S, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true), dt);
                if (r.S.Speed >= 0.9 * top)
                {
                    return i * dt;
                }
            }
            return DartDouble.Infinity;
        }
        // La montura terrestre más chica y la más grande del Códice.
        var land = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Mount == MountKind.Land).ToList();
        land.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(a.MaxSize, b.MaxSize));
        var small = CreatureGenome.Create(((SpeciesDef)(object)land.First), 1L);
        var big = CreatureGenome.Create(((SpeciesDef)(object)land.Last), 1L);
        Comprobar.Test("arranca con peso: nada de 0 a tope al instante; la grande tarda más", () =>
        {
            double ts = timeToSprint(small);
            double tb = timeToSprint(big);
            Comprobar.Expect(ts, Comprobar.GreaterThan(0.5));
            Comprobar.Expect(tb, Comprobar.GreaterThan(ts));
            Comprobar.Expect(tb, Comprobar.LessThan(3L));
        });
        Comprobar.Test("a toda carrera, un giro de 180° traza una curva (no pivota)", () =>
        {
            foreach (var g in DartList<CreatureGenome>.Of(new CreatureGenome[] { small, big }))
            {
                (FlightPhysics P, FlightState S) r = rider(g);
                for (long i = 0; i < 600; i++)
                {
                    r.P.Step(r.S, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true), dt);
                }
                double maxRate = 0.0;
                var last = r.S.Forward.Clone();
                for (long i = 0; i < 600; i++)
                {
                    r.P.Step(r.S, new FlightInput(walk: Vector3.Create(-1.0, 0.0, 0.0), boost: true), dt);
                    var f = r.S.Forward;
                    double a = System.Math.Acos(D.Clamp((double)f.Dot(last), -1.0, 1.0)) / dt;
                    // Aceleración de lado = giro × rapidez, con el tope del agarre.
                    maxRate = System.Math.Max(maxRate, a * System.Math.Abs(r.S.Speed));
                    last = f.Clone();
                }
                Comprobar.Expect(maxRate, Comprobar.LessThanOrEqualTo(MountTuning.Grip(g) * 1.01));
                Comprobar.Expect(r.S.Forward.X, Comprobar.LessThan(-0.95), reason: "terminó dada vuelta");
            }
        });
        Comprobar.Test("la esquiva montada es lateral: no cambia hacia dónde mira", () =>
        {
            (FlightPhysics P, FlightState S) r = rider(small);
            for (long i = 0; i < 240; i++)
            {
                r.P.Step(r.S, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0)), dt);
            }
            var f0 = r.S.Forward.Clone();
            var p0 = r.S.Position.Clone();
            r.P.Step(r.S, new FlightInput(walk: Vector3.Create(0.0, 0.0, 1.0), dodge: true), dt);
            for (long i = 0; i < 60; i++)
            {
                r.P.Step(r.S, new FlightInput(), dt);
            }
            Comprobar.Expect(r.S.Forward.Dot(f0), Comprobar.GreaterThan(0.99));
            var moved = r.S.Position - p0;
            var side = r.S.Up.Cross(f0);
            Comprobar.Expect(System.Math.Abs(moved.Dot(side)), Comprobar.GreaterThan(0.5));
        });
    }
}
