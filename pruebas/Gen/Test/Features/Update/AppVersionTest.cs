// Traducido de test/features/update/app_version_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Update;

public static partial class AppVersionTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la versión del juego es la que lleva el .exe", () =>
        {
            var preset = new DartFile("export_presets.cfg").ReadAsStringSync();
            var m = new DartRegExp("^application/product_version=\"([^\"]+)\\.0\"", multiLine: true).FirstMatch(preset);
            Comprobar.Expect(m, Comprobar.IsNotNull);
            Comprobar.Expect(AppVersionLib.AppVersion, m.Group(1L), reason: "Exporta con tools/exportar.sh, que cambia las dos");
            Comprobar.Expect(SemVer.TryParse(AppVersionLib.AppVersion), Comprobar.IsNotNull);
        });
    }
}
