// Traducido de test/features/combat/surrender_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class SurrenderTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la cansada cae en tres tiempos (§18.13)", () =>
        {
            Comprobar.Expect(Surrender.StageAt(0.0), SurrenderStage.Reel);
            Comprobar.Expect(Surrender.StageAt(0.34), SurrenderStage.Reel);
            Comprobar.Expect(Surrender.StageAt(0.5), SurrenderStage.Sink);
            Comprobar.Expect(Surrender.StageAt(1.0), SurrenderStage.Down);
            Comprobar.Expect(Surrender.StageAt(30.0), SurrenderStage.Down);
            Comprobar.Expect(Surrender.FinalSlowScale, Comprobar.LessThan(0.5));
        });
        Comprobar.Test("gastada bajo el 30 %: más lenta, cabeza baja, resopla más", () =>
        {
            Comprobar.Expect(Surrender.Worn(1.0), 0L);
            Comprobar.Expect(Surrender.Worn(0.3), 0L);
            Comprobar.Expect(Surrender.Worn(0.15), Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(Surrender.Worn(0.0), 1L);
            Comprobar.Expect(Surrender.SpeedScale(0.0), 1L);
            Comprobar.Expect(Surrender.SpeedScale(1.0), Comprobar.CloseTo(0.75, 1e-9));
            Comprobar.Expect(Surrender.BreathEvery(1.0), Comprobar.LessThan(Surrender.BreathEvery(0.0)));
            Comprobar.Expect(Surrender.HeadDrop(1.0), Comprobar.GreaterThan(Surrender.HeadDrop(0.2)));
        });
    }
}
