// Traducido de test/features/update/app_version_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Update;

public static partial class AppVersionTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("app_version.dart coincide con la línea version: del pubspec", () =>
        {
            var pubspec = new DartFile("pubspec.yaml").ReadAsStringSync();
            var m = new DartRegExp("^version:\\s*([^\\s+]+)", multiLine: true).FirstMatch(pubspec);
            Comprobar.Expect(m, Comprobar.IsNotNull);
            Comprobar.Expect(AppVersionLib.AppVersion, m.Group(1L), reason: "Corre tool/release.ps1 (o actualiza lib/app/app_version.dart)");
            Comprobar.Expect(SemVer.TryParse(AppVersionLib.AppVersion), Comprobar.IsNotNull);
        });
    }
}
