// Traducido de test/features/creatures/companion_flight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CompanionFlightTestLib
{

    // Las alas se usan (`criaturas.md` §17.13.1).
    public static void MainOf()
    {
        CompanionLift why(double dist = 3.0, double playerAlt = 0.0, bool water = false, double gap = 0.0, bool stretching = false)
        {
            return CompanionFlight.Why(dist: dist, playerAlt: playerAlt, goalOverWater: water, heightGap: gap, stretching: stretching);
        }
        Comprobar.Test("el Cachorro alado vuela; las que se montan, todavía no", () =>
        {
            var pup = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Name == "Cachorro alado");
            Comprobar.Expect(CompanionFlight.Flies(pup), Comprobar.IsTrue);
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                // (La que se monta por su cuerpo ya volaba a tu lado: sigue.)
                if (s.Rideable && (!s.MountByBody))
                {
                    Comprobar.Expect(CompanionFlight.Flies(s), Comprobar.IsFalse, reason: s.Name);
                }
                if (!s.Wings)
                {
                    Comprobar.Expect(CompanionFlight.Flies(s), Comprobar.IsFalse, reason: s.Name);
                }
            }
        });
        Comprobar.Test("despega por lejos, agua, desnivel o contigo en el aire", () =>
        {
            Comprobar.Expect(why(), CompanionLift.None);
            Comprobar.Expect(why(dist: 20.0), CompanionLift.CatchUp);
            Comprobar.Expect(why(water: true), CompanionLift.Water);
            Comprobar.Expect(why(gap: -4.0), CompanionLift.Drop);
            Comprobar.Expect(why(playerAlt: 10.0), CompanionLift.WithYou);
            Comprobar.Expect(why(stretching: true), CompanionLift.Stretch);
        });
        Comprobar.Test("ya en el aire, te alcanza del todo antes de aterrizar", () =>
        {
            CompanionLift flying(double dist)
            {
                return CompanionFlight.Why(dist: dist, playerAlt: 0.0, goalOverWater: false, heightGap: 0.0, stretching: false, flying: true);
            }
            Comprobar.Expect(flying(10.0), CompanionLift.CatchUp);
            Comprobar.Expect(flying(3.0), CompanionLift.None);
        });
        Comprobar.Test("contigo en el aire vuela a tu altura; sin motivo, aterriza", () =>
        {
            Comprobar.Expect(CompanionFlight.GoalHeight(CompanionLift.WithYou, 20.0), 19.5);
            Comprobar.Expect(CompanionFlight.GoalHeight(CompanionLift.None, 20.0), 0L);
            Comprobar.Expect(CompanionFlight.GoalHeight(CompanionLift.WithYou, 0.0), Comprobar.GreaterThan(CreatureFlight.TakeOff));
            Comprobar.Expect(CompanionFlight.GoalHeight(CompanionLift.Stretch, 0.0), Comprobar.GreaterThan(CreatureFlight.TakeOff));
        });
        Comprobar.Test("te alcanza aunque vayas rápido montado", () =>
        {
            Comprobar.Expect(CompanionFlight.Speed(0.5, 20.0, 10.0), Comprobar.GreaterThan(20L));
            Comprobar.Expect(CompanionFlight.Speed(0.5, 0.0, 0.5), Comprobar.LessThan(5L));
        });
        Comprobar.Test("vuelos cortos de vez en cuando, no seguido", () =>
        {
            Comprobar.Expect(CompanionFlight.NextStretch(0.0), Comprobar.GreaterThanOrEqualTo(20L));
            Comprobar.Expect(CompanionFlight.NextStretch(1.0), Comprobar.LessThanOrEqualTo(70L));
        });
    }
}
