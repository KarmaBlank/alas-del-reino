// Traducido de test/features/flight/stick_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;

public static partial class StickTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la zona muerta quita la deriva y no salta", () =>
        {
            Comprobar.Expect(StickLib.StickDeadzone(0.1, 0.1), (0.0, 0.0));
            var (x, y) = StickLib.StickDeadzone(0.2, 0.0);
            Comprobar.Expect(x, Comprobar.CloseTo(0.0244, 0.001));
            Comprobar.Expect(y, 0L);
            var (fx, _) = StickLib.StickDeadzone(1.0, 0.0);
            Comprobar.Expect(fx, Comprobar.CloseTo(1L, 1e-9));
            // En diagonal a fondo no pasa de 1.
            var (dx, dy) = StickLib.StickDeadzone(1.0, 1.0);
            Comprobar.Expect(dx * dx + dy * dy, Comprobar.CloseTo(1L, 1e-9));
        });
    }
}
