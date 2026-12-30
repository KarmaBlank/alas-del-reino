// Traducido de test/features/update/semver_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Update;

public static partial class SemverTestLib
{

    public static void MainOf()
    {
        SemVer v(string s)
        {
            return SemVer.TryParse(s);
        }
        Comprobar.Test("parsea con y sin v, prerelease y build", () =>
        {
            Comprobar.Expect(v("v1.2.3").ToString(), "1.2.3");
            Comprobar.Expect(v("1.2.3").ToString(), "1.2.3");
            Comprobar.Expect(v(" V0.10.0 ").ToString(), "0.10.0");
            Comprobar.Expect(v("1.0.0-beta.2").Prerelease, DartList<string>.Of(new string[] { "beta", "2" }));
            Comprobar.Expect(v("1.0.0+7"), v("1.0.0"));
            Comprobar.Expect(v("1.0.0-rc.1+abc").ToString(), "1.0.0-rc.1");
        });
        Comprobar.Test("basura → null, sin lanzar", () =>
        {
            foreach (var s in DartList<string>.Of(new string[]
            {
                null,
                "",
                "v",
                "latest",
                "1.2",
                "1.2.3.4",
                "v1.2.x",
                "01.2.3",
                "1.2.3-",
                "v1.2.3 beta",
                "nightly-2026",
                "-1.0.0",
            }))
            {
                Comprobar.Expect(SemVer.TryParse(s), Comprobar.IsNull, reason: $"{D.S(s)}");
            }
        });
        Comprobar.Test("orden numérico (no alfabético)", () =>
        {
            Comprobar.Expect(v("0.10.0") > v("0.9.9"), Comprobar.IsTrue);
            Comprobar.Expect(v("1.0.0") > v("0.99.99"), Comprobar.IsTrue);
            Comprobar.Expect(v("0.1.1") > v("0.1.0"), Comprobar.IsTrue);
            Comprobar.Expect(v("0.1.0") > v("0.1.0"), Comprobar.IsFalse);
            Comprobar.Expect(v("0.1.0").CompareTo(v("v0.1.0")), 0L);
        });
        Comprobar.Test("prerelease: menor que la final y orden SemVer", () =>
        {
            var ordered = DartList<string>.Of(new string[]
            {
                "1.0.0-alpha",
                "1.0.0-alpha.1",
                "1.0.0-alpha.beta",
                "1.0.0-beta",
                "1.0.0-beta.2",
                "1.0.0-beta.11",
                "1.0.0-rc.1",
                "1.0.0",
            }).Map(v).ToList();
            for (long i = 0; i + 1 < ordered.Length; i++)
            {
                Comprobar.Expect(ordered[i] < ordered[i + 1], Comprobar.IsTrue, reason: $"{D.S(ordered[i])} < {D.S(ordered[i + 1])}");
            }
            Comprobar.Expect(v("1.0.0-rc.1") > v("0.9.0"), Comprobar.IsTrue);
        });
    }
}
