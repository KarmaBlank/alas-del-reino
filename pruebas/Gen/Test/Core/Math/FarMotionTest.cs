// Traducido de test/core/math/far_motion_test.dart.
#nullable disable
namespace Worldloom.Test.Core.Math;

public static partial class FarMotionTestLib
{

    /// <summary>
    /// Lo lejano se redibuja antes de moverse un quinto de píxel en 4K
    /// (`rendimiento.md` §10.19).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("entre dos dibujos nunca avanza más de 0,2 píxeles", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 1.0, 50.0, 300.0, 3000.0 }))
            {
                foreach (double v in DartList<double>.Of(new double[] { 0.5, 1.5, 8.0 }))
                {
                    Comprobar.Expect(((FarMotion.Period(d, v) * v) / d) * 2000L, Comprobar.CloseTo(0.2, 1e-9));
                }
            }
        });
        Comprobar.Test("al lado, en cada cuadro; quieto o comparando, sin espera", () =>
        {
            Comprobar.Expect(FarMotion.Period(0.0, 1.0), 0L);
            Comprobar.Expect(FarMotion.Period(500.0, 0.0), 0L);
            FarMotion.Always = true;
            Comprobar.AddTearDown(() => FarMotion.Always = false);
            Comprobar.Expect(FarMotion.Period(3000.0, 1.0), 0L);
        });
    }
}
