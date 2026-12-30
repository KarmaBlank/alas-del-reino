// Traducido de test/features/player/roll_pose_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class RollPoseTestLib
{

    /// <summary>La voltereta hecha bolita (`flight.md` «Momentum a pie»).</summary>
    public static void MainOf()
    {
        Comprobar.Test("empieza de pie y termina de pie, en vueltas enteras", () =>
        {
            foreach (long turns in DartList<long>.Of(new long[] { RollPose.TumbleTurns, RollPose.DodgeTurns }))
            {
                Comprobar.Expect(RollPose.Spin(0.0, turns), Comprobar.CloseTo(0L, 1e-12));
                Comprobar.Expect(RollPose.Spin(1.0, turns), Comprobar.CloseTo(2L * System.Math.PI * turns, 1e-9));
            }
        });
        Comprobar.Test("gira continuo hacia adelante: despacio al empezar, rápido en medio", () =>
        {
            double last = -1.0;
            for (long i = 0; i <= 100; i++)
            {
                double a = RollPose.Spin((double)i / 100, 2L);
                Comprobar.Expect(a, Comprobar.GreaterThan(last));
                last = a;
            }
            double rate(double u)
            {
                return (RollPose.Spin(u + 0.01, 2L) - RollPose.Spin(u, 2L)) / 0.01;
            }
            Comprobar.Expect(rate(0.5), Comprobar.GreaterThan(rate(0.0) * 3L));
        });
        Comprobar.Test("la bolita rueda casi sin patinar en la esquiva de ~2 u", () =>
        {
            double rolled = 2L * System.Math.PI * RollPose.Radius * RollPose.DodgeTurns;
            Comprobar.Expect(rolled, Comprobar.InInclusiveRange(1.6, 2.6));
        });
        Comprobar.Test("la coronilla no se hunde: cabe en la bolita", () =>
        {
            // Del centro de la bolita al cuello (0,098 del modelo) y de ahí a la
            // coronilla (0,054), ya con el mentón al pecho que la acerca.
            const double toNeck = 0.053000000000000005;
            const double head = 0.054;
            double reach = System.Math.Sqrt(toNeck * toNeck + RollPose.CenterFwd * RollPose.CenterFwd) + head * System.Math.Cos(RollPose.Chin * 0.5);
            Comprobar.Expect(reach * TravelerBody.Scale, Comprobar.LessThanOrEqualTo(RollPose.Radius + 0.01));
        });
    }
}
