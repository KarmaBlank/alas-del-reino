// Traducido de test/features/sky/day_cycle_hour_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class DayCycleHourTestLib
{

    public static void MainOf()
    {
        var cycle = new DayCycle();
        var place = cycle.SunDirection(1000.0);
        Comprobar.Test("al mediodía local el sol pasa justo arriba", () =>
        {
            Comprobar.Expect(cycle.LocalHour(place, 1000.0), Comprobar.CloseTo(12L, 1e-6));
            Comprobar.Expect(cycle.SunDirection(1000.0).Dot(place), Comprobar.CloseTo(1L, 1e-6));
        });
        Comprobar.Test("pedir una hora da esa hora, moviendo el reloj lo mínimo", () =>
        {
            foreach (double h in DartList<double>.Of(new double[] { 0.0, 6.5, 17.3, 23.9 }))
            {
                double t = cycle.SecondsForLocalHour(place, 1000.0, h);
                Comprobar.Expect(cycle.LocalHour(place, t), Comprobar.CloseTo(h, 1e-6));
                Comprobar.Expect(System.Math.Abs((t - 1000L)), Comprobar.LessThanOrEqualTo((cycle.DayLength / 2L) + 1e-6));
            }
        });
        Comprobar.Test("a las 18 el sol está en el horizonte", () =>
        {
            double t = cycle.SecondsForLocalHour(place, 1000.0, 18.0);
            Comprobar.Expect(cycle.SunDirection(t).Dot(place), Comprobar.CloseTo(0L, 1e-6));
        });
    }
}
