// Traducido de test/features/creatures/flight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class FlightTestLib
{

    /// <summary>`combate.md` §18.19: las salvajes con alas pelean en el aire.</summary>
    public static void MainOf()
    {
        Comprobar.Test("vuelan las de alas; las demás no", () =>
        {
            var grifo = CreatureFamilyLib.SpeciesByNumber(70L);
            var leon = CreatureFamilyLib.SpeciesByNumber(134L);
            Comprobar.Expect(CreatureFlight.CanFly(grifo), Comprobar.IsTrue);
            Comprobar.Expect(CreatureFlight.CanFly(leon), Comprobar.IsTrue);
            // La serpiente emplumada también (`criaturas.md` §17.13: toda ala
            // sirve; antes tenía alas y no volaba).
            Comprobar.Expect(CreatureFlight.CanFly(CreatureFamilyLib.SpeciesByNumber(49L)), Comprobar.IsTrue);
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (!s.Wings)
                {
                    Comprobar.Expect(CreatureFlight.CanFly(s), Comprobar.IsFalse, reason: s.Name);
                }
            }
        });
        Comprobar.Test("despega con la meta alta y aterriza recién cerca del suelo", () =>
        {
            bool f(double g, double b, bool was)
            {
                return CreatureFlight.Airborne(goalAlt: g, bodyAlt: b, was: was);
            }
            Comprobar.Expect(f(1.0, 0.0, false), Comprobar.IsFalse);
            Comprobar.Expect(f(2.0, 0.0, false), Comprobar.IsTrue);
            // Volando, la meta baja pero ella sigue alta: no cae de golpe.
            Comprobar.Expect(f(0.2, 4.0, true), Comprobar.IsTrue);
            Comprobar.Expect(f(0.2, 0.5, true), Comprobar.IsFalse);
            // Sin parpadeo: entre aterrizar y despegar sigue como estaba.
            Comprobar.Expect(f(1.0, 2.0, true), Comprobar.IsTrue);
        });
        Comprobar.Test("en el aire alcanza al ave planeando, no a la picada", () =>
        {
            foreach (double size in DartList<double>.Of(new double[] { 0.5, 1.0, 1.5, 2.5 }))
            {
                double v = CreatureFlight.Speed(size);
                Comprobar.Expect(v, Comprobar.InInclusiveRange(10.0, 15.0));
            }
        });
        Comprobar.Test("la voladora de práctica es un grifo o un león alado territorial", () =>
        {
            var s = SpawnTable.PracticeFlier();
            Comprobar.Expect(CreatureFlight.CanFly(s), Comprobar.IsTrue);
            Comprobar.Expect(s.Plan, BodyPlan.Quadruped);
            Comprobar.Expect(s.Temperament, Temperament.Territorial);
        });
        Comprobar.Test("el cuerpo sube, se mantiene entero y baja a pisar", () =>
        {
            var body = new CreatureBody(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(70L), 3L), ground: new LocalGround());
            body.Airborne = true;
            // 3 s subiendo y avanzando.
            for (long i = 0; i < 180; i++)
            {
                body.DesiredVelocity.SetValues(4.0, 3.0, 0.0);
                body.Step((double)1L / 60L);
            }
            Comprobar.Expect(body.Center.Y, Comprobar.GreaterThan(5L));
            foreach (double v in body.Frames)
            {
                Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue);
            }
            // El lomo va parejo detrás de la cabeza (no cuelga la cola).
            double head = body.Spine.Point(0L).Y;
            double tail = body.Spine.Point(body.Spine.Count - 1).Y;
            Comprobar.Expect(System.Math.Abs((head - tail)), Comprobar.LessThan(body.Genome.Size * 1.2));
            // Las patas recogidas: lejos del suelo.
            foreach (var f in body.Feet)
            {
                Comprobar.Expect(f.Position.Y, Comprobar.GreaterThan(2L));
            }
            // Baja planeando y al tocar fondo deja de volar.
            for (long i = 0; i < 600 && body.Airborne; i++)
            {
                body.DesiredVelocity.SetValues(2.0, -3.0, 0.0);
                body.Step((double)1L / 60L);
                double alt = body.Center.Y;
                if (alt < CreatureFlight.LandBody)
                {
                    body.Airborne = false;
                }
            }
            Comprobar.Expect(body.Airborne, Comprobar.IsFalse);
            for (long i = 0; i < 120; i++)
            {
                body.DesiredVelocity.SetZero();
                body.Step((double)1L / 60L);
            }
            // Ya en el suelo, nada se hunde.
            Comprobar.Expect(body.Center.Y, Comprobar.InInclusiveRange(0.0, 2.0));
            foreach (double v in body.Frames)
            {
                Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue);
            }
        });
    }
}
