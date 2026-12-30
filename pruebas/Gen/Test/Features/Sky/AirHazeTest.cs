// Traducido de test/features/sky/air_haze_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class AirHazeTestLib
{

    public static void MainOf()
    {
        const double fov = 1.0471975511965976;
        const double deg = 0.017453292519943295;
        Comprobar.Test("a ras de suelo mirando el horizonte no cambia", () =>
        {
            foreach (double e in DartList<double>.Of(new double[] { -30.0, -10.0, 0.0, 10.0, 15.0 }))
            {
                Comprobar.Expect(AirHaze.Factor(2.0, e * deg, fov), 1.0, reason: $"elevación {D.S(e)}°");
                Comprobar.Expect(AirHaze.Factor(19.0, e * deg, fov), 1.0, reason: $"elevación {D.S(e)}°");
            }
        });
        Comprobar.Test("mirando arriba desde el suelo se aclara", () =>
        {
            double f = AirHaze.Factor(2.0, 45L * deg, fov);
            Comprobar.Expect(f, Comprobar.CloseTo(0.45, 0.03));
            Comprobar.Expect(AirHaze.Factor(2.0, 80L * deg, fov), Comprobar.LessThan(f));
        });
        Comprobar.Test("en lo alto se aclara y mirando abajo vuelve, sin pasar de 1", () =>
        {
            double front = AirHaze.Factor(400.0, 0.0, fov);
            Comprobar.Expect(front, Comprobar.CloseTo(0.16, 0.03));
            double down = AirHaze.Factor(400.0, (-60L) * deg, fov);
            Comprobar.Expect(down, Comprobar.GreaterThan(front));
            Comprobar.Expect(down, Comprobar.LessThanOrEqualTo(1.0));
            Comprobar.Expect(AirHaze.Factor(3000.0, 80L * deg, fov), AirHaze.Floor);
        });
    }
}
