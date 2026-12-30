// Traducido de test/features/liquid/wet_patch_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;

public static partial class WetPatchTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la tierra mojada crece, sigue oscura con agua encima y se seca", () =>
        {
            var p = new WetPatch(10.0);
            Comprobar.Expect(p.Radius(10.0), WetPatch.StartRadius);
            Comprobar.Expect(p.Radius(10L + WetPatch.GrowTime), Comprobar.CloseTo(WetPatch.FullRadius, 1e-9));
            Comprobar.Expect(p.Radius(11.0), Comprobar.GreaterThan(p.Radius(10.5)));
            // Entra con fundido (nada aparece de golpe).
            Comprobar.Expect(p.Alpha(10.0), 0L);
            p.WetAt = 10.2;
            Comprobar.Expect(p.Alpha(10.2), Comprobar.CloseTo(WetPatch.Darkness, 1e-9));
            // Mientras el charco sigue ahí, no se aclara.
            p.WetAt = 18.0;
            Comprobar.Expect(p.Alpha(18.0), Comprobar.CloseTo(WetPatch.Darkness, 1e-9));
            // Después se aclara de a poco y se va.
            Comprobar.Expect(p.Alpha(18L + (WetPatch.DryTime / 2L)), Comprobar.InExclusiveRange(0L, WetPatch.Darkness));
            Comprobar.Expect(p.Done(18L + 5.0), Comprobar.IsFalse);
            Comprobar.Expect(p.Done(18L + WetPatch.DryTime), Comprobar.IsTrue);
        });
    }
}
